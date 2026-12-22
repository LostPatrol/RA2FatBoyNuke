#pragma once
#include "Commandlets/Commandlet.h"
#include "NukeAuthor.generated.h"

UCLASS()
class UNukeAuthorCommandlet : public UCommandlet
{
    GENERATED_BODY()
public:
    int32 Main(const FString& Params) override;
};
